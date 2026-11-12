using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media.Imaging;
using Clipboard = System.Windows.Clipboard;

namespace SecureClipboard.Services;

/// <summary>
/// Reads/writes the Windows clipboard with retries — the clipboard
/// can be briefly locked by whichever app last wrote to it.
/// </summary>
public static class ClipboardIo
{
    public static string? ReadText() =>
        Retry(() => Clipboard.ContainsText() ? Clipboard.GetText() : null);

    public static byte[]? ReadImagePng()
    {
        var img = Retry<BitmapSource?>(() =>
            Clipboard.ContainsImage() ? Clipboard.GetImage() : null);
        return img == null ? null : ImageUtil.EncodePng(img);
    }

    public static void WriteText(string text) =>
        RetryVoid(() => Clipboard.SetText(text));

    public static void WriteImage(byte[] png) =>
        RetryVoid(() => Clipboard.SetImage(ImageUtil.Decode(png)));

    private static T? Retry<T>(Func<T?> action)
    {
        for (var i = 0; i < 5; i++)
        {
            try { return action(); }
            catch (ExternalException) { Thread.Sleep(40); }
        }
        return default;
    }

    private static void RetryVoid(Action action)
    {
        for (var i = 0; i < 5; i++)
        {
            try { action(); return; }
            catch (ExternalException) { Thread.Sleep(40); }
        }
    }
}
