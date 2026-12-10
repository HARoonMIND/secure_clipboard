using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows;
using SecureClipboard.Native;
using SecureClipboard.Services;
using WinForms = System.Windows.Forms;

namespace SecureClipboard;

public partial class App : System.Windows.Application
{
    private Mutex? _mutex;
    private MessageWindow? _msg;
    private ClipboardHistory? _history;
    private MainWindow? _popup;
    private WinForms.NotifyIcon? _tray;
    private AppSettings _settings = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        if (e.Args.Contains("--uninstall"))
        {
            ShortcutService.Uninstall();
            Shutdown();
            return;
        }

        _mutex = new Mutex(true, @"Local\SecureClipboard.SingleInstance", out var created);
        if (!created)
        {
            Shutdown();
            return;
        }

        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _settings = SettingsService.Load();
        ThemeManager.Mode = _settings.Theme;
        ThemeManager.Apply();

        _history = new ClipboardHistory(new StorageService())
        {
            MaxItems = _settings.MaxItems
        };
        _history.Load();

        _msg = new MessageWindow();
        _msg.ClipboardUpdated += OnClipboardUpdated;
        _msg.HotkeyPressed += () => _popup!.TogglePopup();
        if (!_msg.RegisterHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey))
            System.Windows.MessageBox.Show(
                $"Could not register the hotkey {_settings.HotkeyDisplay} — " +
                "another app may be using it. Change it in Settings.",
                "Secure Clipboard", MessageBoxButton.OK, MessageBoxImage.Warning);

        _popup = new MainWindow(_history, _msg, OpenSettings, ToggleTheme);
        _history.SuggestionDetected += _ => _tray?.ShowBalloonTip(5000,
            "Secure Clipboard",
            "Password-like text was copied — click to save it securely",
            WinForms.ToolTipIcon.Info);
        CreateTrayIcon();

        // Portable mode: make sure there's a Start-menu icon and an
        // Uninstall entry in Settings → Apps. MSIX handles its own.
        if (!NativeMethods.IsPackaged && !ShortcutService.StartMenuLinkExists)
        {
            try { ShortcutService.Install(); } catch { }
        }

        base.OnStartup(e);
    }

    private void OnClipboardUpdated()
    {
        try
        {
            var text = ClipboardIo.ReadText();
            if (!string.IsNullOrEmpty(text))
            {
                _history!.AddText(text);
                return;
            }
            if (ClipboardIo.ReadImagePng() is { } png)
                _history!.AddImage(png);
        }
        catch { }
    }

    private void OpenSettings()
    {
        var dlg = new SettingsWindow(_settings);
        if (dlg.ShowDialog() != true) return;

        _settings = dlg.Result;
        SettingsService.Save(_settings);
        SettingsService.ApplyStartup(_settings.RunAtStartup);
        ThemeManager.Mode = _settings.Theme;
        ThemeManager.Apply();
        _popup!.UpdateThemeIcon();
        _history!.MaxItems = _settings.MaxItems;
        _history.TrimExcess();
        _history.Save();

        if (!_msg!.RegisterHotkey(_settings.HotkeyModifiers, _settings.HotkeyKey))
            System.Windows.MessageBox.Show(
                $"Could not register {_settings.HotkeyDisplay} — it may be in use by another app.",
                "Secure Clipboard", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void ToggleTheme()
    {
        _settings.Theme = ThemeManager.Toggle();
        SettingsService.Save(_settings);
    }

    private void CreateTrayIcon()
    {
        _tray = new WinForms.NotifyIcon
        {
            Text = "Secure Clipboard",
            Icon = Icon.ExtractAssociatedIcon(Environment.ProcessPath!)
                   ?? CreateLockIcon(),
            Visible = true
        };

        var menu = new WinForms.ContextMenuStrip();
        menu.Items.Add($"Open ({_settings.HotkeyDisplay})", null,
            (_, _) => _popup!.TogglePopup());
        menu.Items.Add("Settings…", null, (_, _) => OpenSettings());
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add("Clear history", null,
            (_, _) => _history!.ClearNonPinned());
        menu.Items.Add("Exit", null, (_, _) => Shutdown());
        _tray.ContextMenuStrip = menu;
        _tray.DoubleClick += (_, _) => _popup!.TogglePopup();
        _tray.BalloonTipClicked += (_, _) =>
        {
            if (_popup!.IsVisible) _popup.Hide();
            else _popup.TogglePopup();
        };
    }

    private static Icon CreateLockIcon()
    {
        var bmp = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var color = Color.FromArgb(0x4C, 0x8D, 0xFF);
            using var pen = new Pen(color, 4);
            using var brush = new SolidBrush(color);
            // shackle
            g.DrawArc(pen, 10, 3, 12, 14, 180, 180);
            // body
            g.FillRectangle(brush, 8, 14, 16, 13);
            // keyhole
            using var hole = new SolidBrush(Color.FromArgb(0x1E, 0x1E, 0x28));
            g.FillEllipse(hole, 14, 18, 4, 4);
        }
        return Icon.FromHandle(bmp.GetHicon());
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        _msg?.Dispose();
        _mutex?.ReleaseMutex();
        base.OnExit(e);
    }
}
