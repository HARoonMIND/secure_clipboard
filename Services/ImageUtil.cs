using System.IO;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace SecureClipboard.Services;

public static class ImageUtil
{
    /// <summary>Decodes PNG bytes into a frozen BitmapSource.</summary>
    public static BitmapSource Decode(byte[] png, int decodeWidth = 0)
    {
        var bi = new BitmapImage();
        bi.BeginInit();
        bi.CacheOption = BitmapCacheOption.OnLoad;
        if (decodeWidth > 0) bi.DecodePixelWidth = decodeWidth;
        bi.StreamSource = new MemoryStream(png);
        bi.EndInit();
        bi.Freeze();
        return bi;
    }

    public static byte[] EncodePng(BitmapSource source)
    {
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(source));
        using var ms = new MemoryStream();
        enc.Save(ms);
        return ms.ToArray();
    }

    public static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data));
}
