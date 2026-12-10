using System.Diagnostics;
using System.IO;
using Microsoft.Win32;
using SecureClipboard.Native;

namespace SecureClipboard.Services;

/// <summary>
/// Portable-mode shell integration: a Start-menu shortcut plus an
/// "Uninstall" entry under Settings → Apps → Installed apps. Everything
/// lives under HKCU so no admin rights are needed. Unused when running
/// as an MSIX package — Windows manages shortcuts/removal there.
/// </summary>
public static class ShortcutService
{
    private const string UninstallKeyPath =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\SecureClipboard";

    public static string StartMenuLinkPath { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
        "Programs", "Secure Clipboard.lnk");

    public static bool StartMenuLinkExists => File.Exists(StartMenuLinkPath);

    /// <summary>
    /// Creates the Start-menu shortcut and registers the app under
    /// Installed apps so Windows offers a normal Uninstall action.
    /// </summary>
    public static void Install()
    {
        var exe = Environment.ProcessPath!;

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StartMenuLinkPath)!);
            var shell = (dynamic)Activator.CreateInstance(
                Type.GetTypeFromProgID("WScript.Shell")!)!;
            var shortcut = shell.CreateShortcut(StartMenuLinkPath);
            shortcut.TargetPath = exe;
            shortcut.WorkingDirectory = AppContext.BaseDirectory;
            shortcut.IconLocation = exe;
            shortcut.Description =
                "Clipboard history with a locked, encrypted secure section";
            shortcut.Save();
        }
        catch { }

        using var key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath);
        key.SetValue("DisplayName", "Secure Clipboard");
        key.SetValue("DisplayIcon", $"\"{exe}\"");
        key.SetValue("InstallLocation", AppContext.BaseDirectory.TrimEnd('\\'));
        key.SetValue("Publisher", "HARoonMIND");
        key.SetValue("DisplayVersion", "1.0.0");
        key.SetValue("UninstallString", $"\"{exe}\" --uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    /// <summary>Removes registry entries, shortcuts, app data and the exe.</summary>
    public static void Uninstall()
    {
        try { Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false); } catch { }
        SettingsService.ApplyStartup(false);
        foreach (var p in Process.GetProcessesByName("SecureClipboard"))
            if (p.Id != Environment.ProcessId)
            {
                try { p.Kill(); } catch { }
            }

        // A running exe can't delete itself — finish the filesystem
        // cleanup from a detached cmd once this process has exited.
        var exe = Environment.ProcessPath!;
        var cmdline = "/c timeout /t 2 /nobreak >nul"
            + $" & del /f /q \"{StartMenuLinkPath}\""
            + $" & rmdir /s /q \"{StorageService.RootDir}\""
            + $" & del /f /q \"{exe}\"";
        Process.Start(new ProcessStartInfo("cmd.exe", cmdline)
            { CreateNoWindow = true, UseShellExecute = false });
    }
}
