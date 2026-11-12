using System.Windows;
using System.Windows.Media;
using Microsoft.Win32;
using MediaColor = System.Windows.Media.Color;

namespace SecureClipboard.Services;

/// <summary>
/// Applies the Light/Dark palette by swapping brush resources on
/// Application.Current.Resources. Windows bind via DynamicResource,
/// so all open windows re-theme immediately.
/// </summary>
public static class ThemeManager
{
    /// <summary>"System", "Light" or "Dark".</summary>
    public static string Mode = "System";

    public static bool IsLight => Mode switch
    {
        "Light" => true,
        "Dark" => false,
        _ => SystemIsLight()
    };

    /// <summary>Reads the Windows "apps use light theme" personalization setting.</summary>
    public static bool SystemIsLight()
    {
        try
        {
            var v = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1);
            return v is int i && i == 1;
        }
        catch { return true; }
    }

    /// <summary>Toggles between explicit Light and Dark. Returns the new mode.</summary>
    public static string Toggle()
    {
        Mode = IsLight ? "Dark" : "Light";
        Apply();
        return Mode;
    }

    /// <summary>Re-resolves and applies the palette (call when Mode changes).</summary>
    public static void Apply()
    {
        var r = System.Windows.Application.Current.Resources;
        var light = IsLight;

        SetBrush(r, "BgWindow",    light ? "#F8FFFFFF" : "#F51E1E28");
        SetBrush(r, "BgCard",      light ? "#FFF0F0F6" : "#FF2A2A3A");
        SetBrush(r, "BgCardHover", light ? "#FFE6E6F0" : "#FF333346");
        SetBrush(r, "BgChip",      light ? "#FFE3E3EC" : "#FF37374A");
        SetBrush(r, "BgChipHover", light ? "#FFD2D2E0" : "#FF4A4A60");
        SetBrush(r, "BgInput",     light ? "#FFF0F0F6" : "#FF2A2A3A");
        SetBrush(r, "FgPrimary",   light ? "#FF1E1E28" : "#FFEAEAF2");
        SetBrush(r, "FgMuted",     light ? "#FF55556A" : "#FF9A9AA5");
        SetBrush(r, "FgDim",       light ? "#FF88889A" : "#FF7D7D90");
        SetBrush(r, "AccentBrush", light ? "#FF2F6FD8" : "#FF4C8DFF");
        SetBrush(r, "OnAccentBrush", "#FFFFFFFF");
        SetBrush(r, "BorderBrush", light ? "#FFD9D9E4" : "#FF3F3F52");
    }

    private static void SetBrush(ResourceDictionary r, string key, string hex) =>
        r[key] = new SolidColorBrush(
            (MediaColor)System.Windows.Media.ColorConverter.ConvertFromString(hex));
}
