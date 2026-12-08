using System.IO;
using System.Text.Json;
using Microsoft.Win32;
using SecureClipboard.Native;

namespace SecureClipboard.Services;

public class AppSettings
{
    public uint HotkeyModifiers { get; set; } =
        NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
    public uint HotkeyKey { get; set; } = 0x56; // V
    public string HotkeyDisplay { get; set; } = "Ctrl+Alt+V";
    public int MaxItems { get; set; } = 30;
    public bool RunAtStartup { get; set; }

    /// <summary>"System", "Light" or "Dark".</summary>
    public string Theme { get; set; } = "System";
}

public static class SettingsService
{
    private const string RunKeyPath =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "SecureClipboard";

    private static readonly string SettingsFile =
        Path.Combine(StorageService.RootDir, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFile))
                return JsonSerializer.Deserialize<AppSettings>(
                    File.ReadAllText(SettingsFile)) ?? new AppSettings();
        }
        catch { }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(StorageService.RootDir);
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(settings));
    }

    /// <summary>Adds/removes the app from the per-user Run key.</summary>
    public static void ApplyStartup(bool enable)
    {
        // Packaged (MSIX) builds autostart via the StartupTask declared in the
        // manifest instead — a Run-key entry would point at the versioned
        // WindowsApps path and break on every update.
        if (NativeMethods.IsPackaged) return;
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
            if (key == null) return;
            if (enable)
                key.SetValue(RunValueName, $"\"{Environment.ProcessPath}\"");
            else
                key.DeleteValue(RunValueName, throwOnMissingValue: false);
        }
        catch { }
    }
}
