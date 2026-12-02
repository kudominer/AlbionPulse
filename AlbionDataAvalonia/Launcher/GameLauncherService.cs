using AlbionDataAvalonia.Settings;
using Avalonia.Threading;
using Microsoft.Win32;
using Serilog;
using System;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace AlbionDataAvalonia.Launcher;

public class GameLauncherService : IDisposable
{
    private readonly SettingsManager _settingsManager;
    private readonly object _timerLock = new();
    private Timer? _processWatcherTimer;
    private int _isPolling;
    private volatile bool _lastGameRunningState;
    private bool _disposed;

    public bool IsGameRunning => _lastGameRunningState;

    public event Action<bool>? GameRunningStateChanged;
    public event Action? GameDetected;

    public GameLauncherService(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
    }

    public void StartProcessWatcher()
    {
        lock (_timerLock)
        {
            if (_disposed || _processWatcherTimer != null)
            {
                return;
            }

            // Poll on a ThreadPool timer so process enumeration never runs on the UI thread.
            _processWatcherTimer = new Timer(_ => PollGameProcess(), null, TimeSpan.Zero, TimeSpan.FromSeconds(3));
        }

        Log.Information("Game process watcher started.");
    }

    public void StopProcessWatcher()
    {
        lock (_timerLock)
        {
            _processWatcherTimer?.Dispose();
            _processWatcherTimer = null;
        }
    }

    private void PollGameProcess()
    {
        if (_disposed || Interlocked.Exchange(ref _isPolling, 1) != 0)
        {
            return;
        }

        try
        {
            var currentRunning = CheckIsGameRunning();

            if (currentRunning != _lastGameRunningState)
            {
                _lastGameRunningState = currentRunning;
                Log.Information("Game running state changed: {IsRunning}", currentRunning);

                Dispatcher.UIThread.Post(() =>
                {
                    GameRunningStateChanged?.Invoke(currentRunning);
                    if (currentRunning)
                    {
                        GameDetected?.Invoke();
                    }
                });
            }
        }
        finally
        {
            Interlocked.Exchange(ref _isPolling, 0);
        }
    }

    public bool CheckIsGameRunning()
    {
        // Compliance: only check process name presence via OS process snapshot;
        // NEVER open handles to read MainModule/memory of Albion Online / BattlEye.
        return HasProcess("Albion-Online")
            || HasProcess("Albion-Online_BE")
            || HasProcess("AlbionLauncher");
    }

    private static bool HasProcess(string processName)
    {
        Process[]? processes = null;
        try
        {
            processes = Process.GetProcessesByName(processName);
            return processes.Length > 0;
        }
        catch (Exception ex)
        {
            Log.Verbose(ex, "Error checking game running process {ProcessName}.", processName);
            return false;
        }
        finally
        {
            if (processes != null)
            {
                foreach (var proc in processes)
                {
                    proc.Dispose();
                }
            }
        }
    }

    public string? DetectGameExecutablePath()
    {
        // 1. Check user configured path first
        if (!string.IsNullOrWhiteSpace(_settingsManager.UserSettings.GameExecutablePath) &&
            File.Exists(_settingsManager.UserSettings.GameExecutablePath))
        {
            return _settingsManager.UserSettings.GameExecutablePath;
        }

        // 2. Common Standalone locations
        string[] commonPaths =
        [
            @"C:\Program Files\AlbionOnline\game\Albion-Online.exe",
            @"C:\Program Files\AlbionOnline\launcher\AlbionLauncher.exe",
            @"C:\Program Files (x86)\AlbionOnline\game\Albion-Online.exe",
            @"C:\Program Files (x86)\AlbionOnline\launcher\AlbionLauncher.exe",
            @"D:\AlbionOnline\game\Albion-Online.exe",
            @"D:\AlbionOnline\launcher\AlbionLauncher.exe",
            @"E:\AlbionOnline\game\Albion-Online.exe",
            @"E:\AlbionOnline\launcher\AlbionLauncher.exe",
        ];

        foreach (var path in commonPaths)
        {
            if (File.Exists(path))
            {
                _settingsManager.UserSettings.GameExecutablePath = path;
                return path;
            }
        }

        // 3. Steam Installation detection
        if (OperatingSystem.IsWindows())
        {
            try
            {
                using var steamKey = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                var steamPath = steamKey?.GetValue("SteamPath") as string;
                if (!string.IsNullOrWhiteSpace(steamPath))
                {
                    var steamGame = Path.Combine(steamPath, "steamapps", "common", "Albion Online", "game", "Albion-Online.exe");
                    if (File.Exists(steamGame))
                    {
                        _settingsManager.UserSettings.GameExecutablePath = steamGame;
                        return steamGame;
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Verbose(ex, "Failed to read Steam registry for Albion Online.");
            }
        }

        return null;
    }

    public bool LaunchGame(out string message)
    {
        if (CheckIsGameRunning())
        {
            message = "Albion Online is already running.";
            return true;
        }

        var exePath = DetectGameExecutablePath();
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
        {
            message = "Could not locate Albion-Online.exe. Please specify game path in Settings.";
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                WorkingDirectory = Path.GetDirectoryName(exePath) ?? string.Empty,
                UseShellExecute = true
            };

            Process.Start(startInfo);
            message = "Albion Online launched successfully!";
            Log.Information("Game launched from {Path}", exePath);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to launch game executable: {Path}", exePath);
            message = $"Failed to launch game: {ex.Message}";
            return false;
        }
    }

    public bool CreateDesktopShortcut(out string message)
    {
        if (!OperatingSystem.IsWindows())
        {
            message = "Desktop shortcut creation is only supported on Windows.";
            return false;
        }

        try
        {
            var desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            var shortcutPath = Path.Combine(desktopDir, "AlbionPulse & Game.lnk");

            var currentExePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(currentExePath))
            {
                using var currentProc = Process.GetCurrentProcess();
                currentExePath = currentProc.MainModule?.FileName;
            }

            if (string.IsNullOrWhiteSpace(currentExePath))
            {
                message = "Could not determine current executable path.";
                return false;
            }

            var escapedShortcut = shortcutPath.Replace("'", "''");
            var escapedExe = currentExePath.Replace("'", "''");
            var escapedWorkDir = (Path.GetDirectoryName(currentExePath) ?? string.Empty).Replace("'", "''");

            var psScript = $"$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut('{escapedShortcut}'); $s.TargetPath = '{escapedExe}'; $s.WorkingDirectory = '{escapedWorkDir}'; $s.IconLocation = '{escapedExe},0'; $s.Description = 'AlbionPulse & Albion Online Assistant'; $s.Save()";

            var startInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{psScript}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            };

            using var proc = Process.Start(startInfo);
            proc?.WaitForExit(5000);

            if (File.Exists(shortcutPath))
            {
                message = "Shortcut 'AlbionPulse & Game' created on Desktop successfully!";
                Log.Information("Desktop shortcut created at {Path}", shortcutPath);
                return true;
            }

            message = "Failed to create desktop shortcut.";
            return false;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to create desktop shortcut");
            message = $"Error: {ex.Message}";
            return false;
        }
    }

    public void Dispose()
    {
        lock (_timerLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _processWatcherTimer?.Dispose();
            _processWatcherTimer = null;
        }
    }
}
