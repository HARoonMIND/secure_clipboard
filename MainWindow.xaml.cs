using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using SecureClipboard.Models;
using SecureClipboard.Native;
using SecureClipboard.Services;
using Button = System.Windows.Controls.Button;
using Brush = System.Windows.Media.Brush;

namespace SecureClipboard;

public partial class MainWindow : Window
{
    private readonly ClipboardHistory _history;
    private readonly MessageWindow _msg;
    private readonly Action _openSettings;
    private readonly Action _toggleTheme;
    private readonly ICollectionView _view;

    private IntPtr _previousForeground;
    private string _tab = "all";
    private bool _sessionVerified;
    private bool _verifying;

    public MainWindow(ClipboardHistory history, MessageWindow msg,
        Action openSettings, Action toggleTheme)
    {
        InitializeComponent();
        _history = history;
        _msg = msg;
        _openSettings = openSettings;
        _toggleTheme = toggleTheme;

        _view = CollectionViewSource.GetDefaultView(_history.Items);
        _view.SortDescriptions.Add(new SortDescription(nameof(ClipItem.IsPinned), ListSortDirection.Descending));
        _view.SortDescriptions.Add(new SortDescription(nameof(ClipItem.Timestamp), ListSortDirection.Descending));
        _view.Filter = FilterItem;
        ClipList.ItemsSource = _view;
        _history.SuggestionDetected += _ => UpdateSuggestionBanner();
        UpdateThemeIcon();
    }

    public void UpdateThemeIcon() =>
        ThemeButton.Content = ThemeManager.IsLight ? "☀" : "☾";

    // ---------- show / hide ----------

    public void TogglePopup()
    {
        if (IsVisible) { HidePopup(); return; }

        // Re-resolve the palette so System mode tracks OS theme changes.
        if (ThemeManager.Mode == "System") ThemeManager.Apply();
        UpdateThemeIcon();

        _previousForeground = NativeMethods.GetForegroundWindow();
        SearchBox.Text = "";
        SetTab("all");
        _view.Refresh();
        UpdateEmptyState();
        UpdateSuggestionBanner();

        PositionAtCursor();
        Show();
        Activate();
        ClipList.SelectedIndex = _view.IsEmpty ? -1 : 0;
        Keyboard.Focus(SearchBox);
    }

    private void HidePopup()
    {
        Hide();
        _sessionVerified = false;
        foreach (var item in _history.Items)
            item.IsRevealed = false;
    }

    /// <summary>
    /// Windows Hello / PIN check — asked once per popup session,
    /// then cached until the popup closes.
    /// </summary>
    private async Task<bool> EnsureVerified()
    {
        if (_sessionVerified) return true;
        if (_verifying) return false; // a prompt is already up
        _verifying = true;
        try
        {
            _sessionVerified = await WindowsHello.VerifyAsync(
                "Verify it's you to access Secure Clipboard secrets");
            return _sessionVerified;
        }
        finally { _verifying = false; }
    }

    private void PositionAtCursor()
    {
        // Position in physical pixels so it lands right under the mouse
        // even on scaled displays.
        var handle = new WindowInteropHelper(this).EnsureHandle();
        var dpi = VisualTreeHelper.GetDpi(this);
        int w = (int)(Width * dpi.DpiScaleX), h = (int)(Height * dpi.DpiScaleY);

        NativeMethods.GetCursorPos(out var p);
        var wa = System.Windows.Forms.Screen
            .FromPoint(new System.Drawing.Point(p.X, p.Y)).WorkingArea;

        int x = p.X - w / 2, y = p.Y + 14;
        x = Math.Clamp(x, wa.Left, Math.Max(wa.Left, wa.Right - w));
        y = y + h > wa.Bottom ? p.Y - h - 14 : y;
        y = Math.Clamp(y, wa.Top, Math.Max(wa.Top, wa.Bottom - h));

        NativeMethods.SetWindowPos(handle, NativeMethods.HWND_TOPMOST,
            x, y, 0, 0, NativeMethods.SWP_NOSIZE);
    }

    // ---------- filtering ----------

    private bool FilterItem(object obj)
    {
        var item = (ClipItem)obj;
        if (_tab == "secure" && !item.IsSecret) return false;
        var q = SearchBox?.Text?.Trim();
        if (!string.IsNullOrEmpty(q))
        {
            if (!item.IsText) return false;
            if (!item.Text.Contains(q, StringComparison.OrdinalIgnoreCase)) return false;
        }
        return true;
    }

    private void SetTab(string tab)
    {
        _tab = tab;
        var accent = (Brush)FindResource("AccentBrush");
        var chip = (Brush)FindResource("BgChip");
        var onAccent = (Brush)FindResource("OnAccentBrush");
        var fg = (Brush)FindResource("FgPrimary");
        TabAll.Background = tab == "all" ? accent : chip;
        TabAll.Foreground = tab == "all" ? onAccent : fg;
        TabSecure.Background = tab == "secure" ? accent : chip;
        TabSecure.Foreground = tab == "secure" ? onAccent : fg;
    }

    private void UpdateEmptyState() =>
        EmptyText.Visibility = _view.IsEmpty ? Visibility.Visible : Visibility.Collapsed;

    private void UpdateSuggestionBanner()
    {
        var s = _history.Suggested;
        SuggestBanner.Visibility =
            s != null && !s.IsSecret && _history.Items.Contains(s)
                ? Visibility.Visible : Visibility.Collapsed;
    }

    private void SuggestLock_Click(object sender, RoutedEventArgs e)
    {
        if (_history.Suggested is { } item) _history.ToggleSecret(item);
        UpdateSuggestionBanner();
        e.Handled = true;
    }

    private void SuggestDismiss_Click(object sender, RoutedEventArgs e)
    {
        _history.ClearSuggestion();
        UpdateSuggestionBanner();
        e.Handled = true;
    }

    // ---------- paste ----------

    private async void Paste(ClipItem item)
    {
        if (item.IsSecret && !await EnsureVerified()) return;
        try
        {
            _msg.IgnoreNextClipboardUpdate();
            if (item.IsText) ClipboardIo.WriteText(item.Text);
            else if (_history.GetImageBytes(item) is { } png) ClipboardIo.WriteImage(png);
            else return;
        }
        catch { return; }

        var target = _previousForeground;
        var own = new WindowInteropHelper(this).Handle;
        HidePopup();

        if (target != IntPtr.Zero && target != own)
        {
            NativeMethods.SetForegroundWindow(target);
            await Task.Delay(120);
            NativeMethods.SendCtrlV();
        }
    }

    // ---------- event handlers ----------

    private void ClipList_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        // Clicks on item buttons are handled by the buttons themselves.
        if (FindAncestor<Button>(e.OriginalSource as DependencyObject) != null) return;
        var lbi = FindAncestor<ListBoxItem>(e.OriginalSource as DependencyObject);
        if (lbi?.DataContext is ClipItem item) Paste(item);
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                HidePopup();
                e.Handled = true;
                break;
            case Key.Enter:
                if (ClipList.SelectedItem is ClipItem sel) Paste(sel);
                e.Handled = true;
                break;
            case Key.Delete:
                if (ClipList.SelectedItem is ClipItem del) _history.Remove(del);
                e.Handled = true;
                break;
        }
    }

    private void SearchBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Down && ClipList.Items.Count > 0)
        {
            ClipList.SelectedIndex = Math.Max(0, ClipList.SelectedIndex);
            ClipList.Focus();
            if (ClipList.ItemContainerGenerator.ContainerFromIndex(ClipList.SelectedIndex)
                is ListBoxItem lbi)
                lbi.Focus();
            e.Handled = true;
        }
        else if (e.Key == Key.Enter && !_view.IsEmpty)
        {
            if (_view.CurrentItem is ClipItem item) Paste(item);
            e.Handled = true;
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _view?.Refresh();
        UpdateEmptyState();
    }

    private void TabAll_Click(object sender, RoutedEventArgs e)
    {
        SetTab("all");
        _view.Refresh();
        UpdateEmptyState();
    }

    private void TabSecure_Click(object sender, RoutedEventArgs e)
    {
        SetTab("secure");
        _view.Refresh();
        UpdateEmptyState();
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        _history.ClearNonPinned();
        UpdateEmptyState();
    }

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        _openSettings();
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        _toggleTheme();
        UpdateThemeIcon();
    }

    private async void Reveal_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } item)
        {
            // Only verification when revealing — hiding again is free.
            if (!item.IsRevealed && !await EnsureVerified()) { e.Handled = true; return; }
            item.IsRevealed = !item.IsRevealed;
        }
        e.Handled = true;
    }

    private async void Lock_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } item)
        {
            // Turning a secret back into a plain item exposes it — verify.
            if (item.IsSecret && !await EnsureVerified()) { e.Handled = true; return; }
            _history.ToggleSecret(item);
        }
        e.Handled = true;
    }

    private void Pin_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } item)
        {
            _history.TogglePin(item);
            _view.Refresh();
        }
        e.Handled = true;
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (ItemOf(sender) is { } item) _history.Remove(item);
        e.Handled = true;
    }

    private void Window_Deactivated(object sender, EventArgs e)
    {
        // Don't collapse while the Windows Hello prompt has focus.
        if (Environment.GetEnvironmentVariable("SC_DEMO") == null
            && IsVisible && !_verifying) HidePopup();
    }

    // ---------- helpers ----------

    private static ClipItem? ItemOf(object sender) =>
        (sender as FrameworkElement)?.DataContext as ClipItem;

    private static T? FindAncestor<T>(DependencyObject? d) where T : DependencyObject
    {
        while (d != null)
        {
            if (d is T t) return t;
            d = VisualTreeHelper.GetParent(d);
        }
        return null;
    }
}
