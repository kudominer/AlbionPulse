using AlbionDataAvalonia.Settings;
using Microsoft.Win32;
using Serilog;
using System;
using System.Diagnostics;
using System.IO;

namespace AlbionDataAvalonia.Launcher;

/// <summary>
/// Strictly passive-compliant game launcher helper:
/// - ZERO process enumeration, ZERO process watchers, ZERO handles opened to game/BattlEye processes.
/// - Always resolves and launches the official Albion Online Launcher (AlbionLauncher.exe) so BattlEye
///   initializes cleanly and never rejects the session for bypassing the launcher.
/// </summary>
public class GameLauncherService
{
    private readonly SettingsManager _settingsManager;

    public GameLauncherService(SettingsManager settingsManager)
    {
        _settingsManager = settingsManager;
    }

    /// <summary>
    /// Returns true if the given path points directly to the game client or BattlEye wrapper
    /// instead of the official AlbionLauncher.exe.
    /// </summary>
    public static bool IsDirectGameClientPath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        var fileName = Path.GetFileName(path.Trim());
        return string.Equals(fileName, "Albion-Online.exe", StringComparison.OrdinalIgnoreCase)
            || string.Equals(fileName, "Albion-Online_BE.exe", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Automatically migrates an existing UserSettings.GameExecutablePath that pointed directly
    /// to game\Albion-Online.exe (or Albion-Online_BE.exe) to the sibling launcher\AlbionLauncher.exe.
    /// </summary>
    public bool NormalizeConfiguredLauncherPath()
    {
        var current = _settingsManager.UserSettings.GameExecutablePath;
        if (!IsDirectGameClientPath(current))
        {
            return false;
        }

        var resolved = TryFindSiblingOfficialLauncher(current) ?? FindInstalledOfficialLauncher();
        if (string.IsNullOrWhiteSpace(resolved) || !File.Exists(resolved))
        {
            return false;
        }

        _settingsManager.UserSettings.GameExecutablePath = resolved;
        Log.Information("Normalized game executable path from direct client to official launcher: {Path}", resolved);
        return true;
    }

    public string? DetectGameExecutablePath()
    {
        // 1. Respect configured path if it already points to a valid non-direct launcher executable
        var configured = _settingsManager.UserSettings.GameExecutablePath;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            if (IsDirectGameClientPath(configured))
            {
                var siblingLauncher = TryFindSiblingOfficialLauncher(configured);
                if (!string.IsNullOrWhiteSpace(siblingLauncher))
                {
                    _settingsManager.UserSettings.GameExecutablePath = siblingLauncher;
                    return siblingLauncher;
                }
            }
            else if (File.Exists(configured))
            {
                return configured;
            }
        }

        // 2. Auto-detect official AlbionLauncher.exe (Standalone / Steam)
        var detected = FindInstalledOfficialLauncher();
        if (!string.IsNullOrWhiteSpace(detected))
        {
            _settingsManager.UserSettings.GameExecutablePath = detected;
            return detected;
        }

        return null;
    }

    public bool LaunchGame(out string message)
    {
        NormalizeConfiguredLauncherPath();

        var configured = _settingsManager.UserSettings.GameExecutablePath;
        if (IsDirectGameClientPath(configured))
        {
            message = "Không thể mở trực tiếp Albion-Online.exe (BattlEye yêu cầu mở qua AlbionLauncher.exe). Hãy chọn đúng AlbionLauncher.exe trong Cài đặt.";
            Log.Warning("Blocked launching direct game client executable to prevent BattlEye kick: {Path}", configured);
            return false;
        }

        var launcherPath = DetectGameExecutablePath();
        if (string.IsNullOrWhiteSpace(launcherPath) || !File.Exists(launcherPath))
        {
            message = "Không tìm thấy AlbionLauncher.exe. Vui lòng chọn đường dẫn AlbionLauncher.exe trong Cài đặt.";
            return false;
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = launcherPath,
                WorkingDirectory = Path.GetDirectoryName(launcherPath) ?? string.Empty,
                UseShellExecute = true
            };

            Process.Start(startInfo);
            message = "Đã mở Albion Online Launcher chính thức!";
            Log.Information("Official Albion Launcher started from {Path}", launcherPath);
            return true;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to launch Albion Launcher: {Path}", launcherPath);
            message = $"Không thể mở Albion Launcher: {ex.Message}";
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
                message = "Could not determine current executable path.";
                return false;
            }

            var escapedShortcut = shortcutPath.Replace("'", "''");
            var escapedExe = currentExePath.Replace("'", "''");
            var escapedWorkDir = (Path.GetDirectoryName(currentExePath) ?? string.Empty).Replace("'", "''");

            var psScript = $"$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut('{escapedShortcut}'); $s.TargetPath = '{escapedExe}'; $s.WorkingDirectory = '{escapedWorkDir}'; $s.IconLocation = '{escapedExe},0'; $s.Description = 'AlbionPulse Passive Market Assistant'; $s.Save()";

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
                message = "Đã tạo shortcut 'AlbionPulse & Game' ngoài Desktop thành công!";
                Log.Information("Desktop shortcut created at {Path}", shortcutPath);
                return true;
            }

            message = "Không thể tạo shortcut ngoài Desktop.";
            return false;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to create desktop shortcut");
            message = $"Error: {ex.Message}";
            return false;
        }
    }

    private static string? TryFindSiblingOfficialLauncher(string directGameExePath)
    {
        try
        {
            var dir = Path.GetDirectoryName(directGameExePath.Trim());
            if (string.IsNullOrWhiteSpace(dir))
            {
                return null;
            }

            // Case 1: ...\AlbionOnline\Albion-Online_BE.exe -> ...\AlbionOnline\launcher\AlbionLauncher.exe
            var directSubLauncher = Path.Combine(dir, "launcher", "AlbionLauncher.exe");
            if (File.Exists(directSubLauncher))
            {
                return directSubLauncher;
            }

            // Case 2: ...\AlbionOnline\game\Albion-Online.exe -> ...\AlbionOnline\launcher\AlbionLauncher.exe
            var parentDir = Directory.GetParent(dir)?.FullName;
            if (!string.IsNullOrWhiteSpace(parentDir))
            {
                var siblingLauncher = Path.Combine(parentDir, "launcher", "AlbionLauncher.exe");
                if (File.Exists(siblingLauncher))
                {
                    return siblingLauncher;
                }
            }
        }
        catch (Exception ex)
        {
            Log.Verbose(ex, "Failed to resolve sibling AlbionLauncher.exe for {Path}", directGameExePath);
        }

        return null;
    }

    private static string? FindInstalledOfficialLauncher()
    {
        // Standalone installations (official AlbionLauncher.exe ONLY — never direct Albion-Online.exe)
        string[] commonLauncherPaths =
        [
            @"C:\Program Files (x86)\AlbionOnline\launcher\AlbionLauncher.exe",
            @"C:\Program Files\AlbionOnline\launcher\AlbionLauncher.exe",
            @"D:\AlbionOnline\launcher\AlbionLauncher.exe",
            @"E:\AlbionOnline\launcher\AlbionLauncher.exe",
        ];

        foreach (var path in commonLauncherPaths)
        {
            if (File.Exists(path))
            {
                return path;
            }
        }

        // Steam installation detection
        if (OperatingSystem.IsWindows())
        {
            try
            {
                using var steamKey = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                var steamPath = steamKey?.GetValue("SteamPath") as string;
                if (!string.IsNullOrWhiteSpace(steamPath))
                {
                    var steamLauncher = Path.Combine(steamPath, "steamapps", "common", "Albion Online", "launcher", "AlbionLauncher.exe");
                    if (File.Exists(steamLauncher))
                    {
                        return steamLauncher;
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
}
