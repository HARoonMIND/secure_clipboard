Add-Type -AssemblyName System.Drawing
Add-Type @'
using System;
using System.Runtime.InteropServices;
public class W32 {
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  public struct RECT { public int Left, Top, Right, Bottom; }
}
'@
$h = [IntPtr]1250288
[W32]::ShowWindow($h, 8) | Out-Null   # SW_SHOWNA (show without activating)
[W32]::SetWindowPos($h, [IntPtr]::Zero, 0, 0, 0, 0, 0x0001 -bor 0x0010) | Out-Null  # topmost
Start-Sleep -Milliseconds 800
$r = New-Object W32+RECT
[W32]::GetWindowRect($h, [ref]$r) | Out-Null
$w = $r.Right - $r.Left + 60; $hh = $r.Bottom - $r.Top + 60
$bmp = New-Object System.Drawing.Bitmap $w, $hh
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.CopyFromScreen($r.Left - 30, $r.Top - 30, 0, 0, $bmp.Size)
$bmp.Save("D:\workspace\experiments\secure_clipboard\screenshots\forced.png")
$g.Dispose(); $bmp.Dispose()
Write-Host "rect $($r.Left),$($r.Top),$($r.Right),$($r.Bottom)"
Write-Host "saved forced.png"
