using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using SecureClipboard.Native;
using SecureClipboard.Services;
using Brush = System.Windows.Media.Brush;

namespace SecureClipboard;

public partial class SettingsWindow : Window
{
    private uint _capturedMods;
    private uint _capturedKey;
    private string _capturedDisplay = "";
    private string _themeChoice;

    public AppSettings Result { get; private set; }

    public SettingsWindow(AppSettings current)
    {
        InitializeComponent();
        Result = current;
        HotkeyBox.Text = current.HotkeyDisplay;
        StartupBox.IsChecked = current.RunAtStartup;
        if (NativeMethods.IsPackaged)
        {
            StartupBox.IsChecked = true;
            StartupBox.IsEnabled = false;
            StartupBox.Content = "Start with Windows (managed by Windows startup apps)";
        }
        else
        {
            PortablePanel.Visibility = Visibility.Visible;
            UpdateStartMenuButton();
        }
        MaxBox.Text = current.MaxItems.ToString();
        _themeChoice = current.Theme;
        MarkThemeChoice();
    }

    private void ThemeChoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement fe && fe.Tag is string tag)
        {
            _themeChoice = tag;
            MarkThemeChoice();
        }
    }

    private void MarkThemeChoice()
    {
        var accent = (Brush)FindResource("AccentBrush");
        var chip = (Brush)FindResource("BgChip");
        var onAccent = (Brush)FindResource("OnAccentBrush");
        var fg = (Brush)FindResource("FgPrimary");
        ThemeSystem.Background = _themeChoice == "System" ? accent : chip;
        ThemeSystem.Foreground = _themeChoice == "System" ? onAccent : fg;
        ThemeLight.Background = _themeChoice == "Light" ? accent : chip;
        ThemeLight.Foreground = _themeChoice == "Light" ? onAccent : fg;
        ThemeDark.Background = _themeChoice == "Dark" ? accent : chip;
        ThemeDark.Foreground = _themeChoice == "Dark" ? onAccent : fg;
    }

    private void HotkeyBox_GotFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        HotkeyBox.Text = "Press a key combination…";
    }

    private void HotkeyBox_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftShift or Key.RightShift
            or Key.LeftAlt or Key.RightAlt or Key.LWin or Key.RWin)
            return;

        var mods = Keyboard.Modifiers;
        if (mods == ModifierKeys.None)
        {
            HotkeyBox.Text = "Hold Ctrl, Alt, Shift or Win plus a key";
            return;
        }

        uint m = 0;
        var parts = new List<string>();
        if (mods.HasFlag(ModifierKeys.Control)) { m |= NativeMethods.MOD_CONTROL; parts.Add("Ctrl"); }
        if (mods.HasFlag(ModifierKeys.Alt)) { m |= NativeMethods.MOD_ALT; parts.Add("Alt"); }
        if (mods.HasFlag(ModifierKeys.Shift)) { m |= NativeMethods.MOD_SHIFT; parts.Add("Shift"); }
        if (mods.HasFlag(ModifierKeys.Windows)) { m |= NativeMethods.MOD_WIN; parts.Add("Win"); }

        _capturedMods = m;
        _capturedKey = (uint)KeyInterop.VirtualKeyFromKey(key);
        parts.Add(key.ToString());
        _capturedDisplay = string.Join("+", parts);
        HotkeyBox.Text = _capturedDisplay;
    }

    private void UpdateStartMenuButton() =>
        StartMenuBtn.Content = ShortcutService.StartMenuLinkExists
            ? "Start menu shortcut — added" : "Add Start menu shortcut";

    private void StartMenu_Click(object sender, RoutedEventArgs e)
    {
        try { ShortcutService.Install(); } catch { }
        UpdateStartMenuButton();
    }

    private void Uninstall_Click(object sender, RoutedEventArgs e)
    {
        if (System.Windows.MessageBox.Show(this,
            "Remove Secure Clipboard? Its Start-menu shortcut, autostart " +
            "entry and all saved clipboard history will be deleted.",
            "Uninstall Secure Clipboard",
            MessageBoxButton.YesNo, MessageBoxImage.Warning) != System.Windows.MessageBoxResult.Yes)
            return;
        ShortcutService.Uninstall();
        System.Windows.Application.Current.Shutdown();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        Result.Theme = _themeChoice;
        if (_capturedKey != 0)
        {
            Result.HotkeyModifiers = _capturedMods;
            Result.HotkeyKey = _capturedKey;
            Result.HotkeyDisplay = _capturedDisplay;
        }
        if (int.TryParse(MaxBox.Text, out var max) && max >= 5 && max <= 500)
            Result.MaxItems = max;
        Result.RunAtStartup = StartupBox.IsChecked == true;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
