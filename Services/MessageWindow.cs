using System.Windows.Interop;
using SecureClipboard.Native;

namespace SecureClipboard.Services;

/// <summary>
/// Hidden message-only window that receives WM_CLIPBOARDUPDATE
/// (clipboard monitor) and WM_HOTKEY (global hotkey) messages.
/// </summary>
public sealed class MessageWindow : IDisposable
{
    private const int HotkeyId = 0x5CB1;

    private readonly HwndSource _source;
    private bool _ignoreNextClipUpdate;

    public event Action? ClipboardUpdated;
    public event Action? HotkeyPressed;

    public IntPtr Handle => _source.Handle;

    public MessageWindow()
    {
        var p = new HwndSourceParameters("SecureClipboardMessageWindow")
        {
            Width = 0,
            Height = 0,
            WindowStyle = 0,
            ParentWindow = NativeMethods.HWND_MESSAGE
        };
        _source = new HwndSource(p);
        _source.AddHook(WndProc);
        NativeMethods.AddClipboardFormatListener(Handle);
    }

    /// <summary>Skips the next clipboard update (raised by our own write).</summary>
    public void IgnoreNextClipboardUpdate() => _ignoreNextClipUpdate = true;

    public bool RegisterHotkey(uint modifiers, uint key)
    {
        NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        return NativeMethods.RegisterHotKey(Handle, HotkeyId,
            modifiers | NativeMethods.MOD_NOREPEAT, key);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        switch (msg)
        {
            case NativeMethods.WM_CLIPBOARDUPDATE:
                if (_ignoreNextClipUpdate) _ignoreNextClipUpdate = false;
                else ClipboardUpdated?.Invoke();
                break;
            case NativeMethods.WM_HOTKEY:
                HotkeyPressed?.Invoke();
                break;
        }
        return IntPtr.Zero;
    }

    public void Dispose()
    {
        NativeMethods.UnregisterHotKey(Handle, HotkeyId);
        NativeMethods.RemoveClipboardFormatListener(Handle);
        _source.Dispose();
    }
}
