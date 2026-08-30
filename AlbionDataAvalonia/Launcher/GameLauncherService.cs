using AlbionDataAvalonia.Settings;
using Avalonia.Threading;
using Microsoft.Win32;
using Serilog;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace AlbionDataAvalonia.Launcher;

public class GameLauncherService
{
    private readonly SettingsManager _settingsManager;
    private DispatcherTimer? _processWatcherTimer;
    private bool _lastGameRunningState;

    public bool IsGameRunning { get; private set; }

    public event Action<bool>? GameRunningStateChanged;
    public event Action? GameDetected;

    public GameLauncherService(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
    }

    public void StartProcessWatcher()
    {
        if (_processWatcherTimer != null) return;

        _lastGameRunningState = CheckIsGameRunning();
        IsGameRunning = _lastGameRunningState;

        _processWatcherTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3)
        };
        _processWatcherTimer.Tick += (s, e) => PollGameProcess();
        _processWatcherTimer.Start();

        Log.Information("Game process watcher started.");
    }

    private void PollGameProcess()
    {
        var currentRunning = CheckIsGameRunning();

        if (currentRunning != _lastGameRunningState)
        {
            _lastGameRunningState = currentRunning;
            IsGameRunning = currentRunning;

            Log.Information("Game running state changed: {IsRunning}", currentRunning);
            GameRunningStateChanged?.Invoke(currentRunning);

            if (currentRunning)
            {
                GameDetected?.Invoke();
            }
        }
    }

    public bool CheckIsGameRunning()
    {
        try
        {
            var p1 = Process.GetProcessesByName("Albion-Online");
            if (p1.Length > 0)
            {
                // Auto-detect and save path if not already set
                TryCapturePathFromProcess(p1[0]);
                return true;
            }

            var p2 = Process.GetProcessesByName("Albion-Online_BE");
            if (p2.Length > 0)
            {
                TryCapturePathFromProcess(p2[0]);
                return true;
            }

            var p3 = Process.GetProcessesByName("AlbionLauncher");
            if (p3.Length > 0)
            {
                TryCapturePathFromProcess(p3[0]);
                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            Log.Verbose(ex, "Error checking game running processes.");
            return false;
        }
    }

    private void TryCapturePathFromProcess(Process process)
    {
        if (string.IsNullOrWhiteSpace(_settingsManager.UserSettings.GameExecutablePath))
        {
            try
            {
                var filePath = process.MainModule?.FileName;
                if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
                {
                    _settingsManager.UserSettings.GameExecutablePath = filePath;
                    Log.Information("Captured game executable path from running process: {Path}", filePath);
                }
            }
            catch { }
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
                currentExePath = Process.GetCurrentProcess().MainModule?.FileName;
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
}
