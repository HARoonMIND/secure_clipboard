using System.Runtime.InteropServices;
using SecureClipboard.Native;

namespace SecureClipboard.Services;

/// <summary>
/// Encrypts/decrypts data with Windows DPAPI (CryptProtectData),
/// scoped to the current Windows user. No key management needed.
/// </summary>
public static class Dpapi
{
    public static byte[] Protect(byte[] data) => Run(data, protect: true);
    public static byte[] Unprotect(byte[] data) => Run(data, protect: false);

    private static byte[] Run(byte[] data, bool protect)
    {
        var inBlob = new NativeMethods.DATA_BLOB
        {
            cbData = data.Length,
            pbData = Marshal.AllocHGlobal(data.Length)
        };
        var outBlob = new NativeMethods.DATA_BLOB();
        try
        {
            Marshal.Copy(data, 0, inBlob.pbData, data.Length);
            bool ok = protect
                ? NativeMethods.CryptProtectData(ref inBlob, "SecureClipboard", IntPtr.Zero,
                    IntPtr.Zero, IntPtr.Zero, NativeMethods.CRYPTPROTECT_UI_FORBIDDEN, ref outBlob)
                : NativeMethods.CryptUnprotectData(ref inBlob, IntPtr.Zero, IntPtr.Zero,
                    IntPtr.Zero, IntPtr.Zero, NativeMethods.CRYPTPROTECT_UI_FORBIDDEN, ref outBlob);
            if (!ok)
                throw new InvalidOperationException(
                    $"DPAPI operation failed (error {Marshal.GetLastWin32Error()})");
            var result = new byte[outBlob.cbData];
            Marshal.Copy(outBlob.pbData, result, 0, outBlob.cbData);
            return result;
        }
        finally
        {
            if (inBlob.pbData != IntPtr.Zero) Marshal.FreeHGlobal(inBlob.pbData);
            if (outBlob.pbData != IntPtr.Zero) NativeMethods.LocalFree(outBlob.pbData);
        }
    }
}
